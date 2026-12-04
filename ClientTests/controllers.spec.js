describe('CourseController', function () {
    var $httpBackend, $controller, $rootScope, $compile, $window;
    var courses = [{ courseId: 1, courseCode: 'CS101', title: 'Programming', credits: 4 }];

    beforeEach(module('courseApp'));

    beforeEach(inject(function (_$httpBackend_, _$controller_, _$rootScope_, _$compile_, _$window_) {
        $httpBackend = _$httpBackend_;
        $controller = _$controller_;
        $rootScope = _$rootScope_;
        $compile = _$compile_;
        $window = _$window_;
        $window.sessionStorage.clear();
        $httpBackend.whenGET(/views\/.*/).respond(200, '');
    }));

    afterEach(function () { $window.sessionStorage.clear(); });

    function create(role) {
        $window.sessionStorage.setItem('role', role);
        return $controller('CourseController');
    }

    it('shows courses after a successful response', function () {
        $httpBackend.expectGET('api/courses').respond(200, courses);

        var vm = create('Student');
        $httpBackend.flush();

        expect(vm.courses).toEqual(courses);
        expect(vm.error).toBeUndefined();
    });

    it('shows an error when loading fails', function () {
        $httpBackend.expectGET('api/courses').respond(500, { message: 'A database error occurred.' });

        var vm = create('Student');
        $httpBackend.flush();

        expect(vm.error).toBe('A database error occurred.');
        expect(vm.courses).toEqual([]);
    });

    it('creates a course, clears the form and reloads', function () {
        $httpBackend.expectGET('api/courses').respond(200, []);
        var vm = create('Teacher');
        $httpBackend.flush();

        vm.form = { courseCode: 'CS101' };
        $httpBackend.expectPOST('api/courses', { courseCode: 'CS101' }).respond(201, {});
        $httpBackend.expectGET('api/courses').respond(200, courses);
        vm.save();
        $httpBackend.flush();

        expect(vm.form).toEqual({});
        expect(vm.courses.length).toBe(1);
    });

    it('keeps the form and shows the reason when saving fails', function () {
        $httpBackend.expectGET('api/courses').respond(200, []);
        var vm = create('Teacher');
        $httpBackend.flush();

        vm.form = { courseCode: 'CS101' };
        $httpBackend.expectPOST('api/courses').respond(409, { message: 'A course with this code already exists.' });
        vm.save();
        $httpBackend.flush();

        expect(vm.error).toBe('A course with this code already exists.');
        expect(vm.form.courseCode).toBe('CS101');
    });

    it('does not delete when the user cancels the confirmation', function () {
        $httpBackend.expectGET('api/courses').respond(200, courses);
        var vm = create('Teacher');
        $httpBackend.flush();
        spyOn($window, 'confirm').and.returnValue(false);

        vm.remove(courses[0]);

        $httpBackend.verifyNoOutstandingRequest();
    });

    describe('role-based view', function () {
        var template;

        // Load the real courses.html so the test breaks if the page stops hiding controls.
        beforeEach(function () {
            var request = new XMLHttpRequest();
            request.open('GET', '/base/CourseApp.Api/wwwroot/views/courses.html', false);
            request.send();
            template = request.responseText;
        });

        function render(role) {
            $httpBackend.expectGET('api/courses').respond(200, courses);
            var scope = $rootScope.$new();
            scope.vm = create(role);
            var element = $compile('<div>' + template + '</div>')(scope);
            $httpBackend.flush();
            return element[0];
        }

        it('hides add, edit and delete controls from a Student', function () {
            var page = render('Student');

            expect(page.querySelector('#course-form')).toBeNull();
            expect(page.querySelector('button.edit')).toBeNull();
            expect(page.querySelector('button.delete')).toBeNull();
            expect(page.textContent).toContain('CS101');
        });

        it('shows add, edit and delete controls to a Teacher', function () {
            var page = render('Teacher');

            expect(page.querySelector('#course-form')).not.toBeNull();
            expect(page.querySelector('button.edit')).not.toBeNull();
            expect(page.querySelector('button.delete')).not.toBeNull();
        });
    });
});
